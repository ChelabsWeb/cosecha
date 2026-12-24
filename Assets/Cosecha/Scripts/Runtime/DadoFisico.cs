// Los d20 de verdad de la mesa del brujo (ROADMAP §8.24; pedido del 15/12: «un d20 con las 20 caras numeradas, tirado
// con física y visto de arriba»). El número ya no se sortea antes: el dado cae con física en la bandeja y sale la cara
// que queda mirando arriba. Acá va la cuenta pura (forma del dado, cara de arriba) y BandejaDados, que arma los
// choques de la bandeja y tira los dados. CasaVista la usa en la sala y los tests la corren con Physics.Simulate.
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha
{
    public static class DadoFisico
    {
        // Con la cara de arriba a menos de ~10° de la vertical el dado está apoyado. Montado sobre un canto, contra la
        // pared o arriba de otro dado queda bastante más torcido (entre dos caras vecinas hay 41,8°).
        public const float Derecho = 0.985f;
        public static bool Apoyado(float plano) => plano >= Derecho;

        // Un d20 de libro, para cuando no hay modelo (los tests): el centro de cada cara, por número. Las opuestas suman 21.
        public static Vector3[] Canonico(float inradio)
        {
            float f = (1 + Mathf.Sqrt(5)) / 2;
            var v = new List<Vector3>();
            foreach (float a in new[] { -1f, 1f })
                foreach (float b in new[] { -f, f }) { v.Add(new Vector3(0, a, b)); v.Add(new Vector3(a, b, 0)); v.Add(new Vector3(b, 0, a)); }
            // caras: tres vértices a una arista (2) de distancia entre sí
            var n = new List<Vector3>();
            for (int i = 0; i < 12; i++)
                for (int j = i + 1; j < 12; j++)
                    for (int k = j + 1; k < 12; k++)
                        if (Arista(v[i], v[j]) && Arista(v[j], v[k]) && Arista(v[i], v[k])) n.Add((v[i] + v[j] + v[k]).normalized);
            var cara = new Vector3[Brujo.Caras + 1];
            var usada = new bool[n.Count]; int num = 1;
            for (int i = 0; i < n.Count; i++)
            {
                if (usada[i]) continue;
                int op = -1; float peor = 0;
                for (int j = 0; j < n.Count; j++) { float d = Vector3.Dot(n[i], n[j]); if (!usada[j] && d < peor) { peor = d; op = j; } }
                usada[i] = usada[op] = true;
                cara[num] = n[i] * inradio; cara[21 - num] = n[op] * inradio; num++;
            }
            return cara;
        }
        static bool Arista(Vector3 a, Vector3 b) => Mathf.Abs((a - b).magnitude - 2f) < 1e-3f;

        // El número de la cara que mira arriba y qué tan derecha quedó (1 = apoyado de lleno).
        public static int Arriba(Quaternion rot, Vector3[] cara, out float plano)
        {
            int mejor = 0; plano = -2;
            for (int k = 1; k < cara.Length; k++)
            {
                float y = (rot * cara[k].normalized).y;
                if (y > plano) { plano = y; mejor = k; }
            }
            return mejor;
        }

        // El giro más corto que deja apoyada la cara que ya está arriba.
        public static Quaternion Enderezar(Quaternion rot, Vector3[] cara)
        {
            int k = Arriba(rot, cara, out _);
            return Quaternion.FromToRotation(rot * cara[k].normalized, Vector3.up) * rot;
        }

        // Un giro cualquiera, parejo en todas las direcciones.
        public static Quaternion GiroAlAzar(System.Random r)
        {
            double u1 = r.NextDouble(), u2 = r.NextDouble() * 2 * System.Math.PI, u3 = r.NextDouble() * 2 * System.Math.PI;
            double a = System.Math.Sqrt(1 - u1), b = System.Math.Sqrt(u1);
            return new Quaternion((float)(a * System.Math.Sin(u2)), (float)(a * System.Math.Cos(u2)), (float)(b * System.Math.Sin(u3)), (float)(b * System.Math.Cos(u3)));
        }

        // La malla de choque: el sólido que encierran los planos de las caras (cara[k] = centro de la cara k). Sale el
        // icosaedro liso, sin el bisel ni los números en relieve del modelo.
        public static Mesh Malla(Vector3[] cara)
        {
            int n = cara.Length - 1;
            float r = cara[1].magnitude, eps = r * 1e-3f;
            var vs = new List<Vector3>();
            for (int i = 1; i <= n; i++)
                for (int j = i + 1; j <= n; j++)
                    for (int k = j + 1; k <= n; k++)
                    {
                        if (!Cruce(cara[i], cara[j], cara[k], out var p)) continue;
                        bool adentro = true;
                        for (int m = 1; m <= n && adentro; m++) adentro = Vector3.Dot(cara[m].normalized, p) <= cara[m].magnitude + eps;
                        if (!adentro) continue;
                        bool nuevo = true;
                        foreach (var q in vs) if ((q - p).sqrMagnitude < eps * eps * 100) { nuevo = false; break; }
                        if (nuevo) vs.Add(p);
                    }
            var ts = new List<int>();
            var en = new List<int>();
            for (int k = 1; k <= n; k++)
            {
                var nk = cara[k].normalized; en.Clear();
                for (int i = 0; i < vs.Count; i++) if (Mathf.Abs(Vector3.Dot(nk, vs[i]) - cara[k].magnitude) < eps * 10) en.Add(i);
                // abanico alrededor del centro, ordenado para que la normal salga hacia afuera
                Vector3 eje = (vs[en[0]] - cara[k]).normalized, otro = Vector3.Cross(nk, eje);
                en.Sort((a, b) => Angulo(vs[a] - cara[k], eje, otro).CompareTo(Angulo(vs[b] - cara[k], eje, otro)));
                for (int i = 1; i + 1 < en.Count; i++) { ts.Add(en[0]); ts.Add(en[i]); ts.Add(en[i + 1]); }
            }
            var mesh = new Mesh { name = "D20Choque" };
            mesh.SetVertices(vs); mesh.SetTriangles(ts, 0); mesh.RecalculateBounds();
            return mesh;
        }
        static float Angulo(Vector3 d, Vector3 eje, Vector3 otro) => Mathf.Atan2(Vector3.Dot(d, otro), Vector3.Dot(d, eje));

        // El punto donde se cruzan tres planos (cada uno pasa por c y es perpendicular a c).
        static bool Cruce(Vector3 a, Vector3 b, Vector3 c, out Vector3 p)
        {
            Vector3 na = a.normalized, nb = b.normalized, nc = c.normalized;
            float det = Vector3.Dot(na, Vector3.Cross(nb, nc));
            if (Mathf.Abs(det) < 1e-4f) { p = default; return false; }
            p = (a.magnitude * Vector3.Cross(nb, nc) + b.magnitude * Vector3.Cross(nc, na) + c.magnitude * Vector3.Cross(na, nb)) / det;
            return true;
        }
    }

    // El golpe de un dado contra el paño, la pared u otro dado, para el sonido.
    public sealed class DadoGolpe : MonoBehaviour
    {
        public System.Action<float> golpe;
        void OnCollisionEnter(Collision c) => golpe?.Invoke(c.relativeVelocity.magnitude);
    }

    // La bandeja con física: un cajón de choques invisibles sobre el paño (piso, cuatro paredes y tapa, para que ningún
    // dado se escape) y los tres d20 con cuerpo rígido: los dos tuyos y el del brujo. Los dados y el cajón solo chocan
    // entre ellos, así la mesa y lo demás de la sala no estorban.
    public sealed class BandejaDados
    {
        public const int Capa = 2;                  // «Ignore Raycast»: las paredes invisibles no frenan los rayos por defecto
        public const float Techo = 0.45f;           // alto del cajón sobre el paño
        public const float Grosor = 0.12f;          // de las paredes: gruesas para que un dado rápido no las cruce
        public const float Limite = 6f;             // segundos: pasado esto, el dado se acomoda solo sobre la cara que tiene arriba
        public const float Arranque = 0.28f;        // de apretar a que salgan tus dados: lo que tarda la cámara en subir
        public const float Demora = 0.25f;          // el brujo tira un poquito después que vos
        const float VelQuieta = 0.03f, GiroQuieto = 0.4f, Calma = 0.2f, Acomodo = 0.22f;
        // Por debajo de esta velocidad un choque no rebota. Tiene que quedar arriba de lo que la gravedad suma en un paso
        // (0,2 m/s): si no, el dado apoyado sigue dando saltitos y no se duerme nunca.
        const float Rebote = 0.6f, Contacto = 0.003f;
        const int Empujones = 3;

        enum Estado { Guardado, Quieto, Esperando, Rodando, Acomodando }
        sealed class D
        {
            public Transform t; public Rigidbody rb; public Renderer[] rs; public Vector3[] cara; public float inradio, circun;
            public Estado e = Estado.Guardado; public int num, empujones; public float edad, calma, espera, k;
            public Vector3 p0, p1, vel, giro; public Quaternion r0, r1;
        }

        readonly D[] dados;
        readonly Vector3 centro, der, frente;
        readonly Vector2 tam;
        readonly GameObject choques;
        readonly List<Object> propios = new List<Object>();
        System.Random azar = new System.Random();
        float umbral = -1;

        public event System.Action<float> Golpe;
        public int Acomodados { get; private set; }  // cuántas veces un dado no se asentó solo y hubo que acomodarlo

        // bandeja: el centro del paño, con forward hacia el brujo. tam: ancho y fondo por dentro. dados: los dos tuyos y
        // el del brujo. caras[i][k]: el centro de la cara k del dado i, en su espacio y en metros.
        public BandejaDados(Transform bandeja, Vector2 tam, Transform[] dados, Vector3[][] caras)
        {
            this.tam = tam; centro = bandeja.position;
            frente = bandeja.forward; frente.y = 0; frente.Normalize(); der = Vector3.Cross(Vector3.up, frente);

            var pano = Material("Pano", 0.32f, 0.6f); var madera = Material("BordeBandeja", 0.45f, 0.4f); var hueso = Material("Dado", 0.45f, 0.38f);
            choques = new GameObject("BandejaChoques") { layer = Capa };
            choques.transform.SetPositionAndRotation(centro, Quaternion.LookRotation(frente, Vector3.up));
            float g = Grosor, w = tam.x + 2 * g, d = tam.y + 2 * g;
            Caja(new Vector3(0, -g / 2, 0), new Vector3(w, g, d), pano);
            Caja(new Vector3(0, Techo + g / 2, 0), new Vector3(w, g, d), madera);
            foreach (float s in new[] { -1f, 1f })
            {
                Caja(new Vector3(s * (tam.x + g) / 2, Techo / 2, 0), new Vector3(g, Techo, d), madera);
                Caja(new Vector3(0, Techo / 2, s * (tam.y + g) / 2), new Vector3(w, Techo, g), madera);
            }

            this.dados = new D[dados.Length];
            for (int i = 0; i < dados.Length; i++)
            {
                if (!dados[i]) continue;
                var x = new D { t = dados[i], cara = caras[i], inradio = caras[i][1].magnitude, rs = dados[i].GetComponentsInChildren<Renderer>(true) };
                x.circun = x.inradio * 1.2584f;
                var malla = DadoFisico.Malla(x.cara); propios.Add(malla);
                // el choque va en un hijo sin escala: la malla ya está en metros
                var hijo = new GameObject("Choque") { layer = Capa }; hijo.transform.SetParent(x.t, false);
                float esc = x.t.lossyScale.x; hijo.transform.localScale = Vector3.one / (esc > 1e-6f ? esc : 1);
                var mc = hijo.AddComponent<MeshCollider>(); mc.convex = true; mc.sharedMesh = malla; mc.sharedMaterial = hueso; mc.excludeLayers = ~(1 << Capa); mc.contactOffset = Contacto;
                x.rb = x.t.GetComponent<Rigidbody>(); if (!x.rb) x.rb = x.t.gameObject.AddComponent<Rigidbody>();
                x.rb.mass = 0.03f; x.rb.linearDamping = 0.05f; x.rb.angularDamping = 0.15f; x.rb.maxAngularVelocity = 60f;
                if (Application.isPlaying) x.rb.interpolation = RigidbodyInterpolation.Interpolate;
                x.rb.isKinematic = true;
                var golpe = x.t.GetComponent<DadoGolpe>(); if (!golpe) golpe = x.t.gameObject.AddComponent<DadoGolpe>();
                golpe.golpe = v => Golpe?.Invoke(v);
                this.dados[i] = x;
                Guardar(i);
            }
        }

        PhysicsMaterial Material(string nombre, float rebote, float roce)
        {
            var m = new PhysicsMaterial(nombre) { bounciness = rebote, dynamicFriction = roce, staticFriction = roce * 1.15f };
            propios.Add(m); return m;
        }

        void Caja(Vector3 c, Vector3 s, PhysicsMaterial m)
        {
            var b = choques.AddComponent<BoxCollider>(); b.center = c; b.size = s; b.sharedMaterial = m; b.excludeLayers = ~(1 << Capa); b.contactOffset = Contacto;
        }

        public void Destruir()
        {
            if (umbral >= 0) { Physics.bounceThreshold = umbral; umbral = -1; }
            if (choques) Object.DestroyImmediate(choques);
            foreach (var o in propios) if (o) Object.DestroyImmediate(o);
            propios.Clear();
        }

        // ---------- dónde está cada cosa ----------
        // En el paño: x a tu derecha, y para arriba, z hacia el brujo.
        public Vector3 Local(Vector3 p) { p -= centro; return new Vector3(Vector3.Dot(p, der), p.y, Vector3.Dot(p, frente)); }
        public Vector3 Mundo(Vector3 l) => centro + der * l.x + Vector3.up * l.y + frente * l.z;

        D De(int i) => i >= 0 && i < dados.Length ? dados[i] : null;
        public bool Visible(int i) { var d = De(i); return d != null && d.e != Estado.Guardado && d.e != Estado.Esperando; }
        public bool Quieto(int i) { var d = De(i); return d != null && d.e == Estado.Quieto; }
        public int Numero(int i) => De(i)?.num ?? 0;
        public Vector3 Pos(int i) { var d = De(i); return d != null ? d.t.position : centro; }
        public float Inradio => De(0)?.inradio ?? 0.03f;
        public bool Rodando { get { foreach (var d in dados) if (d != null && (d.e == Estado.Esperando || d.e == Estado.Rodando || d.e == Estado.Acomodando)) return true; return false; } }

        // ---------- quietos ----------
        void Ver(D d, bool on) { foreach (var r in d.rs) if (r) r.enabled = on; }

        void Frenar(D d)
        {
            if (!d.rb.isKinematic) { d.rb.linearVelocity = Vector3.zero; d.rb.angularVelocity = Vector3.zero; }
            d.rb.collisionDetectionMode = CollisionDetectionMode.Discrete; d.rb.isKinematic = true;
        }

        void Poner(D d, Vector3 p, Quaternion r) { d.t.SetPositionAndRotation(p, r); d.rb.position = p; d.rb.rotation = r; }

        public void Guardar(int i)
        {
            var d = De(i); if (d == null) return;
            Frenar(d); d.rb.detectCollisions = false; Ver(d, false); d.e = Estado.Guardado;
        }

        // Un dado ya quieto con el número pedido arriba (el arranque y las capturas). lugar: un punto del paño.
        public void Reposar(int i, int num, Vector3 lugar, float giro)
        {
            var d = De(i); if (d == null) return;
            Frenar(d); d.rb.detectCollisions = true; Ver(d, true);
            var l = Local(lugar); l.y = d.inradio;
            num = Mathf.Clamp(num, 1, d.cara.Length - 1);
            Poner(d, Mundo(l), Quaternion.AngleAxis(giro, Vector3.up) * Quaternion.FromToRotation(d.cara[num], Vector3.up));
            d.num = num; d.e = Estado.Quieto;
        }

        // ---------- la tirada ----------
        float Entre(float a, float b) => a + (b - a) * (float)azar.NextDouble();
        Vector3 Direccion() => DadoFisico.GiroAlAzar(azar) * Vector3.up;

        // Se levantan los dados de la tirada anterior, los tuyos salen de tu borde hacia el brujo y el suyo viene de
        // enfrente, un poco después. Con ventaja o desventaja tirás dos.
        public void Tirar(Modo m, System.Random azar = null)
        {
            if (azar != null) this.azar = azar;
            if (umbral < 0) { umbral = Physics.bounceThreshold; Physics.bounceThreshold = Rebote; }
            bool dos = Brujo.Dados(m) == 2;
            Lanzar(0, dos ? -0.1f : 0f, dos ? 0.03f : 0.06f, 1, Arranque);
            if (dos) Lanzar(1, 0.1f, 0.03f, 1, Arranque + 0.05f); else Guardar(1);
            Lanzar(2, 0, 0.12f, -1, Arranque + Demora);
            Physics.SyncTransforms();
        }

        void Lanzar(int i, float x, float suelto, float lado, float espera)
        {
            var d = De(i); if (d == null) return;
            Guardar(i);
            d.p0 = Mundo(new Vector3(x + Entre(-suelto, suelto), Entre(0.14f, 0.2f), -lado * (tam.y / 2 - d.circun - 0.03f)));
            d.r0 = DadoFisico.GiroAlAzar(azar);
            d.vel = frente * (lado * Entre(1.3f, 2.0f)) + der * Entre(-0.35f, 0.35f) + Vector3.up * Entre(0.2f, 0.7f);
            d.giro = Direccion() * Entre(14f, 26f);
            d.espera = espera; d.e = Estado.Esperando;
            if (espera <= 0) Soltar(d);
        }

        void Soltar(D d)
        {
            Ver(d, true); Poner(d, d.p0, d.r0);
            d.rb.isKinematic = false; d.rb.detectCollisions = true; d.rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            d.rb.linearVelocity = d.vel; d.rb.angularVelocity = d.giro; d.rb.WakeUp();
            d.e = Estado.Rodando; d.edad = d.calma = 0; d.empujones = 0;
        }

        // Después de cada paso de la física: suelta al que esperaba, mira quién se quedó quieto y, cuando están todos
        // apoyados, lee los números.
        public void Paso(float dt)
        {
            bool falta = false;
            foreach (var d in dados)
            {
                if (d == null) continue;
                if (d.e == Estado.Esperando) { d.espera -= dt; if (d.espera <= 0) Soltar(d); falta = true; }
                else if (d.e == Estado.Acomodando)
                {
                    d.k += dt / Acomodo; float u = Mathf.Clamp01(d.k); u = u * u * (3 - 2 * u);
                    Poner(d, Vector3.Lerp(d.p0, d.p1, u), Quaternion.Slerp(d.r0, d.r1, u));
                    if (d.k >= 1) d.e = Estado.Quieto;
                }
                else if (d.e == Estado.Rodando)
                {
                    d.edad += dt;
                    bool lento = d.rb.linearVelocity.sqrMagnitude < VelQuieta * VelQuieta && d.rb.angularVelocity.sqrMagnitude < GiroQuieto * GiroQuieto;
                    d.calma = lento ? d.calma + dt : 0;
                    var l = Local(d.rb.position);
                    bool afuera = Mathf.Abs(l.x) > tam.x / 2 + 0.01f || Mathf.Abs(l.z) > tam.y / 2 + 0.01f || l.y < -0.01f || l.y > Techo + 0.01f;
                    if (afuera || d.edad > Limite) Acomodar(d);
                }
            }
            bool todos = !falta;
            foreach (var d in dados)
            {
                if (d == null || d.e != Estado.Rodando) continue;
                if (d.calma < Calma) { todos = false; continue; }
                if (BienApoyado(d)) continue;
                todos = false;
                if (d.empujones < Empujones) Empujar(d); else Acomodar(d);
            }
            if (todos)
                foreach (var d in dados)
                    if (d != null && d.e == Estado.Rodando) { d.num = DadoFisico.Arriba(d.rb.rotation, d.cara, out _); Frenar(d); d.e = Estado.Quieto; }
            if (umbral >= 0 && !Rodando) { Physics.bounceThreshold = umbral; umbral = -1; }
        }

        // Sobre una cara y en el paño (no arriba de otro dado).
        bool BienApoyado(D d)
        {
            DadoFisico.Arriba(d.rb.rotation, d.cara, out float plano);
            return DadoFisico.Apoyado(plano) && Mathf.Abs(Local(d.rb.position).y - d.inradio) < 0.004f;
        }

        // Quedó montado en un canto, contra la pared o sobre otro dado: un golpecito para que termine de caer.
        void Empujar(D d)
        {
            d.empujones++; d.calma = 0; d.rb.WakeUp();
            var alCentro = centro - d.rb.position; alCentro.y = 0;
            d.rb.AddForce(Vector3.up * 1.1f + alCentro.normalized * 0.5f, ForceMode.VelocityChange);
            d.rb.AddTorque(Direccion() * 8f, ForceMode.VelocityChange);
        }

        // No se asentó solo: gira lo que falta hasta apoyar la cara que ya tiene arriba, adentro del paño y sin pisar a otro.
        void Acomodar(D d)
        {
            Acomodados++;
            d.p0 = d.rb.position; d.r0 = d.rb.rotation;
            Frenar(d);
            d.num = DadoFisico.Arriba(d.r0, d.cara, out _);
            d.r1 = DadoFisico.Enderezar(d.r0, d.cara);
            var l = Local(d.p0); float mx = tam.x / 2 - d.circun, mz = tam.y / 2 - d.circun;
            for (int vuelta = 0; vuelta < 4; vuelta++)
            {
                l.x = Mathf.Clamp(l.x, -mx, mx); l.z = Mathf.Clamp(l.z, -mz, mz);
                foreach (var o in dados)
                {
                    if (o == null || o == d || o.e == Estado.Guardado || o.e == Estado.Esperando) continue;
                    var lo = Local(o.e == Estado.Acomodando ? o.p1 : o.rb.position);
                    var dif = new Vector2(l.x - lo.x, l.z - lo.z); float min = (d.circun + o.circun) * 1.02f;
                    if (dif.magnitude >= min) continue;
                    if (dif.sqrMagnitude < 1e-8f) dif = Vector2.right;
                    dif = dif.normalized * min; l.x = lo.x + dif.x; l.z = lo.z + dif.y;
                }
            }
            l.y = d.inradio;
            d.p1 = Mundo(l); d.k = 0; d.e = Estado.Acomodando;
        }
    }
}

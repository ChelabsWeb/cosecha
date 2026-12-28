// Qué hace el cuerpo de cada empleado en cada momento: cosechar, llevar el canasto, volcarlo, el tiro de Curri y el remate y el
// festejo de los demás. Funciones puras: a los t segundos de arrancar, dónde van las manos, los pies, la cadera y el torso. Las
// dibuja CuerpoPeon.cs arriba del clip (quieto, caminar, trotar) y las prueban los tests.
// Las medidas son las de Curri (cadera a 1,02 m, hombros a 1,52); CuerpoPeon las lleva al tamaño de cada uno.
using UnityEngine;

namespace Cosecha
{
    // Un brazo: por ángulos (b, z, t, c, como Peones.Pose) o, con «ik», llevando la palma a un lugar.
    public struct PoseBrazo
    {
        public float usa;                   // cuánto manda sobre el braceo del clip, 0..1
        public float ik;                    // 0 = por ángulos, 1 = la palma va a «mano»
        public float b, z, t, c;
        public Vector3 mano;                // la palma, desde el medio de los hombros (x derecha, y arriba, z adelante)
        public Vector3 codo;                // hacia dónde dobla el codo
        public Vector3 dedos, pulgar;       // hacia dónde apuntan los dedos y el pulgar
        public Vector3 cierra;              // grados por falange: índice, los otros tres y pulgar
        public float quiebre;               // grados que se quiebra la muñeca hacia el pulgar

        public static PoseBrazo Lerp(in PoseBrazo x, in PoseBrazo y, float k)
        {
            var r = new PoseBrazo { usa = Mathf.Lerp(x.usa, y.usa, k), cierra = Vector3.Lerp(x.cierra, y.cierra, k), quiebre = Mathf.Lerp(x.quiebre, y.quiebre, k) };
            // el que todavía no pesa nada no arrastra: el brazo entra derecho en la pose nueva
            var a = x.usa < 0.02f ? y : x; var d = y.usa < 0.02f ? x : y;
            r.ik = Mathf.Lerp(a.ik, d.ik, k);
            var a2 = a.ik < 0.02f ? d : a; var d2 = d.ik < 0.02f ? a : d;
            r.mano = Vector3.Lerp(a2.mano, d2.mano, k); r.codo = Vector3.Slerp(a2.codo, d2.codo, k); r.dedos = Vector3.Slerp(a2.dedos, d2.dedos, k); r.pulgar = Vector3.Slerp(a2.pulgar, d2.pulgar, k);
            var a1 = a.ik > 0.98f ? d : a; var d1 = d.ik > 0.98f ? a : d;
            r.b = Mathf.Lerp(a1.b, d1.b, k); r.z = Mathf.Lerp(a1.z, d1.z, k); r.t = Mathf.Lerp(a1.t, d1.t, k); r.c = Mathf.Lerp(a1.c, d1.c, k);
            return r;
        }
    }

    public struct PosePeon
    {
        public PoseBrazo L, R;
        public float adelante, lado, giro;          // el torso, en grados: se inclina, se ladea (a su derecha) y gira (a su derecha)
        public float cabeza, cabezaLado, cabezaGiro;    // ídem la cabeza: positivo mira abajo
        public Vector3 cadera;                      // cuánto se corre la cadera
        public float pies;                          // 1 = los pies van a pieL y pieR; 0 = los lleva el clip
        public Vector3 pieL, pieR;                  // desde donde pisa parado (x derecha, y arriba, z adelante)
        public float puntaL, puntaR;                // grados que levanta la punta del pie
        public float ojos, cejas, boca;             // párpados cerrados 0..1; cejas arriba 0..1; boca abierta 0..1
        public float vuelco;                        // grados que se vuelca el canasto

        public static PosePeon Lerp(in PosePeon a, in PosePeon b, float k, float kPies) => new PosePeon
        {
            L = PoseBrazo.Lerp(a.L, b.L, k), R = PoseBrazo.Lerp(a.R, b.R, k),
            adelante = Mathf.Lerp(a.adelante, b.adelante, k), lado = Mathf.Lerp(a.lado, b.lado, k), giro = Mathf.Lerp(a.giro, b.giro, k),
            cabeza = Mathf.Lerp(a.cabeza, b.cabeza, k), cabezaLado = Mathf.Lerp(a.cabezaLado, b.cabezaLado, k), cabezaGiro = Mathf.Lerp(a.cabezaGiro, b.cabezaGiro, k),
            cadera = Vector3.Lerp(a.cadera, b.cadera, kPies), pies = Mathf.Lerp(a.pies, b.pies, kPies),
            pieL = Vector3.Lerp(a.pieL, b.pieL, kPies), pieR = Vector3.Lerp(a.pieR, b.pieR, kPies),
            puntaL = Mathf.Lerp(a.puntaL, b.puntaL, kPies), puntaR = Mathf.Lerp(a.puntaR, b.puntaR, kPies),
            ojos = Mathf.Lerp(a.ojos, b.ojos, k), cejas = Mathf.Lerp(a.cejas, b.cejas, k), boca = Mathf.Lerp(a.boca, b.boca, k), vuelco = Mathf.Lerp(a.vuelco, b.vuelco, k),
        };
    }

    // Una curva por puntos (segundo, valor), suave entre uno y otro.
    public sealed class Curva
    {
        readonly float[] p;
        public Curva(params float[] puntos) { p = puntos; }
        public float this[float t]
        {
            get
            {
                if (t <= p[0]) return p[1];
                for (int i = 2; i < p.Length; i += 2)
                    if (t < p[i]) { float u = (t - p[i - 2]) / (p[i] - p[i - 2]); return Mathf.Lerp(p[i - 1], p[i + 1], u * u * (3 - 2 * u)); }
                return p[p.Length - 1];
            }
        }
    }

    public static partial class PosesPeon
    {
        public static readonly Vector3 Suelta = new Vector3(12, 16, 6), Puno = new Vector3(64, 68, 32), Abierta = new Vector3(2, 3, -6), Senala = new Vector3(0, 74, 38), Agarra = new Vector3(26, 30, 14);

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        // Un brazo que lleva la palma a un lugar. lado: -1 izquierdo, +1 derecho; las x van «hacia afuera», así los dos se escriben igual.
        static PoseBrazo Ir(float lado, Vector3 mano, Vector3 codo, Vector3 dedos, Vector3 pulgar, Vector3 cierra)
        {
            Vector3 E(Vector3 v) => new Vector3(v.x * lado, v.y, v.z);
            return new PoseBrazo { usa = 1, ik = 1, mano = E(mano), codo = E(codo).normalized, dedos = E(dedos).normalized, pulgar = E(pulgar).normalized, cierra = cierra };
        }
        // Por ángulos, para los que ya estaban probados así.
        static PoseBrazo Ang(float b, float z, float t, float c, Vector3 cierra) => new PoseBrazo { usa = 1, b = b, z = z, t = t, c = c, cierra = cierra };

        static float S(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }

        // ---------- el canasto ----------
        // Lo lleva con las dos manos, a los costados; el paso lo hamaca. vuelco: grados que lo inclina.
        static void Canasto(ref PosePeon p, float alto, float lejos, float vuelco)
        {
            Quaternion q = Quaternion.AngleAxis(vuelco, Vector3.right);
            for (int l = -1; l <= 1; l += 2)
            {
                var a = Ir(l, V(0.185f, alto, lejos), V(0.9f, -0.7f, -0.3f), q * V(-0.1f, -0.35f, 1f), q * V(0f, 1f, 0.35f), Agarra);
                if (l < 0) p.L = a; else p.R = a;
            }
            p.vuelco = vuelco;
        }

        // paso: la fase del paso, 0..1 (dos pasos).
        public static PosePeon Lleva(float paso)
        {
            var p = new PosePeon { adelante = -5, cabeza = 3 };
            Canasto(ref p, -0.4f + 0.012f * Mathf.Sin(paso * 4 * Mathf.PI), 0.35f, 4f * Mathf.Sin(paso * 2 * Mathf.PI));
            return p;
        }

        // Volcarlo en la boca del pistaccio: lo sube, lo da vuelta y lo baja. Dura 0,7 s; a esa altura cobra.
        static readonly Curva vAlto = new Curva(0, -0.38f, 0.3f, 0.02f, 0.7f, 0.04f), vLejos = new Curva(0, 0.35f, 0.3f, 0.42f, 0.7f, 0.46f), vVuelco = new Curva(0.12f, 0, 0.55f, 118f);
        public static PosePeon Vuelca(float t)
        {
            var p = new PosePeon { adelante = -6 + 16 * S(t / 0.5f), cabeza = 6, cejas = 0.4f, pies = 1, pieL = V(-0.03f, 0, 0.16f), pieR = V(0.04f, 0, -0.12f), cadera = V(0, -0.04f, 0.04f) };
            Canasto(ref p, vAlto[t], vLejos[t], vVuelco[t]);
            return p;
        }

        // ---------- cosechar ----------
        // Con la izquierda sostiene el tallo; la derecha corta un cogollo, lo arranca y vuelve por otro.
        public const float Corte = 0.42f;                       // segundos por cogollo
        public static PosePeon Cosecha(float t)
        {
            float u = Mathf.Repeat(t / Corte, 1f), tira = S(u / 0.45f) * (1 - S((u - 0.6f) / 0.4f));
            int n = Mathf.FloorToInt(t / Corte + 0.5f) % 3;     // cambia de cogollo con la mano abajo
            var p = new PosePeon
            {
                adelante = 11 - 3 * tira, giro = -4 + 10 * tira, cabeza = 8, cabezaGiro = 4 * (n - 1), pies = 1, cadera = V(0, -0.045f - 0.02f * tira, 0.05f),
                pieL = V(-0.05f, 0, 0.13f), pieR = V(0.06f, 0, -0.1f),
            };
            p.L = Ir(-1, V(0.07f, -0.22f, 0.47f), V(1f, -0.8f, -0.2f), V(-0.35f, 0.05f, 1f), V(0f, 1f, 0f), Agarra);
            Vector3 arriba = V(0.03f + 0.05f * (n - 1), -0.04f + 0.08f * (n - 1), 0.5f), abajo = V(0.27f, -0.26f, 0.3f);
            p.R = Ir(1, Vector3.Lerp(arriba, abajo, tira), V(1f, -0.7f, -0.3f), V(-0.3f, 0.1f, 1f), V(-0.35f, 1f, 0f), Vector3.Lerp(Suelta, Puno, S(u / 0.15f) * (1 - S((u - 0.6f) / 0.25f))));
            return p;
        }

        // ---------- el tiro de Curri ----------
        // En suspensión: flexiona, sube con la pelota arriba de la frente y suelta con el brazo estirado (a los 0,42 s). La mano
        // queda quebrada, y cae.
        public const float Suelta3 = 0.42f;
        static readonly Curva tCadera = new Curva(0, 0, 0.14f, -0.17f, 0.42f, 0.2f, 0.62f, 0.02f, 0.72f, -0.07f, 0.9f, 0), tPies = new Curva(0.2f, 0, 0.42f, 0.17f, 0.6f, 0);
        static readonly Curva tManoY = new Curva(0, -0.3f, 0.26f, 0.2f, 0.34f, 0.3f, 0.43f, 0.58f), tManoZ = new Curva(0, 0.32f, 0.26f, 0.2f, 0.43f, 0.24f), tQuiebra = new Curva(0.34f, 0, 0.5f, 1);
        public static PosePeon Tira(float t)
        {
            float q = tQuiebra[t], c = tCadera[t], pie = tPies[t];
            var p = new PosePeon
            {
                pies = 1, cadera = V(0, c, 0), pieL = V(-0.03f, pie, 0.02f), pieR = V(0.03f, pie, 0.1f), puntaL = -160f * pie, puntaR = -160f * pie,
                adelante = 8 * S(t / 0.14f) * (1 - S((t - 0.14f) / 0.2f)) - 3, cabeza = -12 * S(t / 0.3f), cejas = 0.5f,
            };
            p.R = Ir(1, V(0.12f, tManoY[t], tManoZ[t]), V(0.25f, -1f, 0.5f), Vector3.Slerp(V(-0.1f, 0.75f, -0.65f), V(0f, -0.35f, 1f), q), V(-1f, 0.1f, 0f), Vector3.Lerp(Abierta, Suelta, q));
            // la izquierda acompaña al costado de la pelota y se abre al soltar
            p.L = Ir(-1, V(0.05f + 0.13f * q, tManoY[Mathf.Min(t, 0.36f)] + 0.02f, tManoZ[t] + 0.02f), V(0.9f, -0.7f, 0.3f), V(-0.1f, 1f, 0.1f), V(0f, 0.1f, -1f), Abierta);
            return p;
        }

        // «Noche, noche»: los ángulos aprobados (Peones.PoseNoche). Los ojos se cierran cuando las manos ya llegaron.
        public static PosePeon Noche(float t)
        {
            var n = Peones.PoseNoche; float e = S(t / 0.25f);
            return new PosePeon
            {
                L = Ang(n.bL, n.zL, n.tL, n.cL, Abierta), R = Ang(n.bR, n.zR, n.tR, n.cR, Abierta), cabeza = n.hA * e, cabezaLado = n.hZ * e, lado = -4 * e,
                pies = 1, cadera = V(-0.03f * e, -0.02f * e, 0), pieR = V(0.03f, 0, 0.05f), ojos = S((t - 0.16f) / 0.1f), cejas = 0.6f * e,
            };
        }

        // ---------- los festejos ----------
        static PosePeon Salta(float t, float ritmo, float alto)
        {
            float s = Mathf.Abs(Mathf.Sin(t * ritmo)), y = alto * s, baja = 0.07f * (1 - s);
            return new PosePeon { pies = 1, cadera = V(0, y - baja, 0), pieL = V(-0.05f, y * 0.8f, 0), pieR = V(0.05f, y * 0.8f, 0), puntaL = -130 * y, puntaR = -130 * y };
        }

        public static PosePeon Festeja(Golpe g, float t)
        {
            PosePeon p;
            switch (g)
            {
                case Golpe.TiroLibre:                           // los dos índices al cielo
                    p = Salta(t, 3f, 0.03f); p.cabeza = -24; p.adelante = -7; p.ojos = 0; p.cejas = 0.8f;
                    for (int l = -1; l <= 1; l += 2)
                    {
                        var a = Ir(l, V(0.3f, 0.55f + 0.02f * Mathf.Sin(t * 6f), 0.05f), V(1f, 0f, -0.3f), V(0f, 1f, 0f), V(-0.4f, 0f, -1f), Senala);
                        if (l < 0) p.L = a; else p.R = a;
                    }
                    return p;
                case Golpe.Bombazo:                             // el puño, para arriba y para abajo, con todo el cuerpo
                    {
                        float s = 0.5f + 0.5f * Mathf.Sin(t * 13f);
                        p = new PosePeon { pies = 1, cadera = V(0, -0.1f * s, 0.02f), pieL = V(-0.08f, 0, 0.18f), pieR = V(0.08f, 0, -0.14f), adelante = 12 * s - 4, giro = -14, cabeza = -8, cejas = 1, boca = 1 };
                        p.R = Ir(1, V(0.3f, Mathf.Lerp(0.42f, 0.02f, s), 0.3f), V(0.8f, -1f, 0f), V(-0.1f, 1f, 0.15f), V(-0.4f, 0f, -1f), Puno);
                        p.L = Ir(-1, V(0.3f, -0.42f, 0.14f), V(1f, 0.1f, -0.7f), V(-0.4f, -0.4f, 1f), V(-0.3f, 1f, 0.2f), Puno);
                        return p;
                    }
                case Golpe.Volea:                               // el arquero: un brazo apunta, el otro tensa la cuerda y suelta
                    {
                        float u = Mathf.Repeat(t, 1.1f), tensa = S((u - 0.1f) / 0.4f), suelta = S((u - 0.66f) / 0.07f);
                        p = new PosePeon { pies = 1, cadera = V(0.03f, -0.07f, -0.03f), pieL = V(-0.12f, 0, 0.2f), pieR = V(0.1f, 0, -0.2f), giro = 34, lado = 5 * tensa, cabezaGiro = -34, cabeza = -7, cejas = 0.7f, boca = suelta };
                        p.L = Ir(-1, V(0.56f, 0.12f, 0.42f), V(0.3f, -1f, 0f), V(0.75f, 0.1f, 0.6f), V(0f, 1f, 0f), Puno);
                        Vector3 cara = V(-0.02f, 0.1f, 0.28f), atras = V(0.27f, 0.12f, 0.1f), ido = V(0.46f, 0.24f, -0.06f);
                        p.R = Ir(1, Vector3.Lerp(Vector3.Lerp(cara, atras, tensa), ido, suelta), V(1f, 0.15f, -0.7f), Vector3.Slerp(V(-1f, 0.05f, 0.45f), V(-0.2f, 1f, 0f), suelta), V(0f, 1f, 0.2f), Vector3.Lerp(Puno, Abierta, suelta));
                        return p;
                    }
                case Golpe.Volcada:                             // saca músculo y ruge
                    {
                        float s = 0.5f + 0.5f * Mathf.Sin(t * 9f);
                        p = new PosePeon { pies = 1, cadera = V(0, -0.12f - 0.02f * s, 0), pieL = V(-0.15f, 0, 0.02f), pieR = V(0.15f, 0, 0.02f), adelante = 6 - 4 * s, cabeza = -10 - 4 * s, cejas = 0, boca = 1 };
                        for (int l = -1; l <= 1; l += 2)
                        {
                            var a = Ir(l, V(0.4f - 0.03f * s, 0.27f + 0.02f * s, 0.05f), V(1f, -0.15f, 0.05f), V(-0.55f, 1f, 0f), V(-0.5f, -0.2f, -1f), Puno);
                            if (l < 0) p.L = a; else p.R = a;
                        }
                        return p;
                    }
                case Golpe.Saque:                               // les abre los brazos a la tribuna
                    p = Salta(t, 2.6f, 0.02f); p.adelante = -10; p.cabeza = -14; p.cabezaGiro = 16 * Mathf.Sin(t * 2.4f); p.cejas = 0.9f;
                    p.L = Ir(-1, V(0.6f, -0.02f, 0.26f), V(0.3f, -1f, -0.3f), V(1f, 0.25f, 0.45f), V(0.3f, 0.1f, -1f), Abierta);
                    p.R = Ir(1, V(0.6f, 0.02f, 0.22f), V(0.3f, -1f, -0.3f), V(0.7f, 0.5f, 0.4f), V(0f, 0.9f, -0.6f), Puno);
                    return p;
                default:                                        // Curri: los dos brazos en V y saltitos
                    p = Salta(t, 7f, 0.1f); p.cabeza = -12; p.cabezaLado = 8 * Mathf.Sin(t * 5f); p.cejas = 0.8f; p.boca = 0.6f;
                    for (int l = -1; l <= 1; l += 2)
                    {
                        var a = Ir(l, V(0.46f, 0.48f + 0.03f * Mathf.Sin(t * 14f), 0.08f), V(1f, -0.5f, 0f), V(0.45f, 1f, 0.05f), V(-0.4f, 0.1f, -1f), Abierta);
                        if (l < 0) p.L = a; else p.R = a;
                    }
                    return p;
            }
        }

        // La erró: las manos a la cabeza.
        public static PosePeon Lamenta(float t)
        {
            float e = S(t / 0.3f);
            var p = new PosePeon { pies = 1, cadera = V(0, -0.1f * e, -0.02f), pieL = V(-0.06f, 0, 0.06f), pieR = V(0.06f, 0, -0.04f), adelante = 14 * e, cabeza = 10 * e, cabezaGiro = 9 * Mathf.Sin(t * 5f) * e, ojos = 0.75f * e, cejas = e, boca = 0.4f * e };
            for (int l = -1; l <= 1; l += 2)
            {
                var a = Ir(l, V(0.15f, 0.33f, 0.04f), V(1f, 0.1f, 0.35f), V(-0.55f, 0.8f, -0.2f), V(0.1f, -0.2f, -1f), Suelta);
                if (l < 0) p.L = a; else p.R = a;
            }
            return p;
        }

        // ---------- los remates ----------
        // La patada, en segundos hasta el golpe (0 = le pega): toma envión para atrás, clava el pie de apoyo al lado de la pelota,
        // la otra pierna va atrás con la rodilla doblada y sale como un látigo.
        static readonly Curva kCadZ = new Curva(-0.7f, 0, -0.42f, -0.34f, 0f, 0.26f, 0.22f, 0.34f), kCadY = new Curva(-0.7f, 0, -0.42f, -0.05f, -0.12f, -0.09f, 0.12f, 0.02f, 0.3f, 0);
        static readonly Curva kApoyoZ = new Curva(-0.6f, 0, -0.4f, -0.42f, -0.34f, -0.42f, -0.12f, 0.44f), kApoyoY = new Curva(-0.6f, 0, -0.5f, 0.09f, -0.4f, 0, -0.34f, 0, -0.23f, 0.13f, -0.12f, 0);
        static readonly Curva kPegaZ = new Curva(-0.7f, 0, -0.5f, -0.4f, -0.3f, -0.42f, -0.1f, -0.42f, 0f, 0.74f, 0.14f, 1f, 0.32f, 0.8f), kPegaY = new Curva(-0.7f, 0, -0.6f, 0.08f, -0.5f, 0, -0.3f, 0, -0.1f, 0.42f, 0f, 0.16f, 0.14f, 0.7f, 0.32f, 0.35f);
        static readonly Curva kTorso = new Curva(-0.7f, 0, -0.35f, 14f, -0.1f, 4f, 0.04f, 15f, 0.25f, 6f), kGiro = new Curva(-0.45f, 0, -0.1f, 22f, 0.08f, -20f, 0.3f, -12f), kPunta = new Curva(-0.3f, 0, -0.1f, -45f, 0f, -38f, 0.2f, -20f);

        // zurda: le pega con la izquierda. fuerza: 1 = tiro libre; más, más abierto y con más torso.
        public static PosePeon Patea(float s, bool zurda, float fuerza)
        {
            float l = zurda ? -1 : 1;                           // el lado de la pierna que pega
            var p = new PosePeon { pies = 1, cadera = V(-0.05f * l, kCadY[s], kCadZ[s]), adelante = kTorso[s] * fuerza, giro = kGiro[s] * l * fuerza, lado = -7 * l * S((s + 0.2f) / 0.2f), cabeza = 22 * (1 - S((s - 0.02f) / 0.2f)), cejas = 0.4f };
            Vector3 pega = V(-0.1f * l * S((s + 0.1f) / 0.1f), kPegaY[s], kPegaZ[s]), apoyo = V(-0.06f * l, kApoyoY[s], kApoyoZ[s]);
            if (zurda) { p.pieL = pega; p.pieR = apoyo; p.puntaL = kPunta[s]; } else { p.pieR = pega; p.pieL = apoyo; p.puntaR = kPunta[s]; }
            // los brazos equilibran: el del lado de apoyo se abre adelante, el otro va atrás; después del golpe se cruzan
            float abre = S((s + 0.4f) / 0.25f), cruza = S((s + 0.02f) / 0.16f);
            var a = Ir(-l, Vector3.Lerp(V(0.32f, -0.45f, 0.1f), Vector3.Lerp(V(0.6f, 0.04f, 0.12f), V(0.4f, -0.12f, 0.34f), cruza), abre), V(0.4f, -0.6f, -1f), V(0.9f, -0.1f, 0.3f), V(0f, 0.5f, 1f), Suelta);
            var b = Ir(l, Vector3.Lerp(V(0.32f, -0.45f, 0.1f), Vector3.Lerp(V(0.5f, -0.2f, 0.16f), V(0.46f, -0.24f, -0.26f), cruza), abre), V(0.5f, -0.2f, -1f), V(0.7f, -0.7f, 0f), V(0f, 0.4f, 1f), Suelta);
            if (zurda) { p.R = a; p.L = b; } else { p.L = a; p.R = b; }
            return p;
        }

        // La volea: la tira para arriba con las dos manos, se echa para atrás y le pega en el aire, a la altura de la cadera.
        static readonly Curva oTira = new Curva(0, -0.38f, 0.12f, -0.46f, 0.26f, 0.12f), oCadZ = new Curva(0.2f, 0, 0.45f, -0.12f, 0.78f, 0.34f, 1.1f, 0.28f), oCadY = new Curva(0, 0, 0.12f, -0.1f, 0.26f, 0, 0.5f, -0.1f, 0.78f, 0.04f, 1.05f, -0.04f);
        static readonly Curva oPegaZ = new Curva(0.3f, 0, 0.55f, -0.42f, 0.66f, -0.38f, 0.78f, 1.2f, 0.92f, 1.05f, 1.08f, 0.55f), oPegaY = new Curva(0.3f, 0, 0.55f, 0.2f, 0.66f, 0.42f, 0.78f, 1.08f, 0.92f, 1.12f, 1.08f, 0.35f);
        static readonly Curva oApoyoZ = new Curva(0.34f, 0, 0.58f, 0.3f), oApoyoY = new Curva(0.34f, 0, 0.46f, 0.1f, 0.58f, 0), oTorso = new Curva(0, 6f, 0.26f, -8f, 0.55f, -4f, 0.78f, -34f, 1.08f, -12f);
        public static PosePeon Volea(float t)
        {
            float abre = S((t - 0.3f) / 0.25f);
            var p = new PosePeon
            {
                pies = 1, cadera = V(-0.05f * abre, oCadY[t], oCadZ[t]), pieR = V(-0.04f, oPegaY[t], oPegaZ[t]), pieL = V(-0.02f, oApoyoY[t], oApoyoZ[t]), puntaR = -40 * S((t - 0.5f) / 0.1f),
                adelante = oTorso[t], giro = 16 * abre * (1 - 2 * S((t - 0.68f) / 0.12f)), lado = -10 * S((t - 0.6f) / 0.18f), cabeza = -16 * S(t / 0.25f) + 14 * S((t - 0.6f) / 0.18f), cejas = 0.6f,
            };
            for (int l = -1; l <= 1; l += 2)
            {
                var a = Ir(l, Vector3.Lerp(V(0.15f, oTira[t], 0.42f), V(0.58f, 0.02f, l < 0 ? 0.18f : -0.12f), abre), V(0.6f, -1f, -0.4f), Vector3.Slerp(V(0f, 0.4f, 1f), V(1f, -0.1f, 0.2f), abre), Vector3.Slerp(V(1f, 0.6f, 0f), V(0f, 0.4f, 1f), abre), Abierta);
                if (l < 0) p.L = a; else p.R = a;
            }
            return p;
        }

        // El saque: la izquierda tira la pelota, flexiona con la raqueta atrás de la espalda y le pega bien arriba (a los 0,52 s).
        static readonly Curva sCadY = new Curva(0, 0, 0.3f, -0.17f, 0.52f, 0.12f, 0.72f, -0.06f), sTorso = new Curva(0, 4f, 0.32f, -20f, 0.52f, 4f, 0.72f, 26f), sPies = new Curva(0.36f, 0, 0.52f, 0.13f, 0.66f, 0);
        static readonly Curva sIzq = new Curva(0, -0.3f, 0.24f, 0.55f, 0.4f, 0.5f, 0.6f, -0.3f);
        public static PosePeon Saque(float t)
        {
            float carga = S((t - 0.05f) / 0.27f), pega = S((t - 0.37f) / 0.15f), baja = S((t - 0.54f) / 0.18f);
            var p = new PosePeon
            {
                pies = 1, cadera = V(0, sCadY[t], 0.06f + 0.12f * pega), pieL = V(-0.02f, sPies[t], 0.2f), pieR = V(0.06f, sPies[t], -0.18f + 0.3f * baja), puntaL = -190 * sPies[t], puntaR = -190 * sPies[t],
                adelante = sTorso[t], giro = 34 * carga * (1 - pega) - 26 * baja, lado = 9 * carga * (1 - pega) - 8 * pega * (1 - baja), cabeza = -28 * carga * (1 - pega) - 14 * pega * (1 - baja), cejas = 0.5f, boca = pega * (1 - baja),
            };
            p.L = Ir(-1, V(0.2f, sIzq[t], Mathf.Lerp(0.3f, 0.16f, carga)), V(0.8f, -0.8f, 0f), Vector3.Slerp(V(0f, 1f, 0.3f), V(0.2f, -0.6f, 1f), pega), V(1f, 0f, -0.2f), Abierta);
            Vector3 abajo = V(0.3f, -0.42f, 0.18f), trofeo = V(0.3f, 0.2f, -0.12f), arriba = V(0.1f, 0.58f, 0.2f), fin = V(-0.2f, -0.36f, 0.4f);
            Vector3 mano = Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(abajo, trofeo, carga), arriba, pega), fin, baja);
            Vector3 dedos = Vector3.Slerp(Vector3.Slerp(Vector3.Slerp(V(0f, -1f, 0.3f), V(-0.2f, 0.75f, -0.55f), carga), V(-0.1f, 1f, 0.12f), pega), V(-0.6f, -0.7f, 0.5f), baja);
            Vector3 pulgar = Vector3.Slerp(Vector3.Slerp(Vector3.Slerp(V(0f, 0.3f, 1f), V(-0.3f, -0.4f, -1f), carga), V(-0.7f, 0.1f, -0.7f), pega), V(-0.5f, 0.2f, -0.6f), baja);
            p.R = Ir(1, mano, V(1f, -0.15f - 0.5f * baja, -0.35f), dedos, pulgar, Puno);
            p.R.quiebre = -44 * pega * (1 - 0.5f * baja);
            return p;
        }

        // La volcada: flexiona, sube con el canasto atrás de la cabeza, lo clava (a los 0,6 s) y se queda colgado hasta el segundo.
        // Lo que sube lo mueve el juego (Peon.alto); acá, el cuerpo.
        static readonly Curva dCad = new Curva(0, 0, 0.18f, -0.3f, 0.32f, 0, 1f, 0, 1.12f, -0.26f, 1.3f, -0.04f), dY = new Curva(0, -0.38f, 0.18f, -0.5f, 0.45f, 0.42f, 0.56f, 0.5f, 0.66f, -0.1f, 1f, -0.04f, 1.15f, -0.4f);
        static readonly Curva dZ = new Curva(0, 0.35f, 0.18f, 0.2f, 0.45f, 0.02f, 0.56f, -0.02f, 0.66f, 0.46f, 1f, 0.42f, 1.15f, 0.25f), dTorso = new Curva(0, 0, 0.18f, 26f, 0.5f, -18f, 0.66f, 34f, 1f, 14f, 1.12f, 20f, 1.3f, 4f);
        static readonly Curva dPieY = new Curva(0.24f, 0, 0.5f, 0.42f, 0.7f, 0.3f, 0.95f, 0.1f, 1.02f, 0), dPieZ = new Curva(0.24f, 0, 0.5f, -0.34f, 0.7f, 0.24f, 0.95f, 0.05f, 1.02f, 0), dVuelco = new Curva(0.2f, 0, 0.5f, -40f, 0.66f, 120f);
        public static PosePeon Volcada(float t)
        {
            var p = new PosePeon
            {
                pies = 1, cadera = V(0, dCad[t], 0), adelante = dTorso[t], pieR = V(0.04f, dPieY[t], dPieZ[t]), pieL = V(-0.04f, 0.55f * dPieY[t], -0.5f * dPieZ[t]), puntaL = -70 * dPieY[t], puntaR = -70 * dPieY[t],
                cabeza = -14 * S((t - 0.2f) / 0.2f) * (1 - S((t - 0.56f) / 0.1f)), boca = S((t - 0.5f) / 0.1f), cejas = 0.2f,
            };
            Canasto(ref p, dY[t], dZ[t], dVuelco[t]);
            return p;
        }

        // El rayo de Bong: un brazo estirado al cielo en diagonal y el otro doblado, los dos índices para el mismo lado.
        public static PosePeon Rayo(float t)
        {
            float late = 0.015f * Mathf.Sin(t * 7f);
            var p = new PosePeon { pies = 1, cadera = V(0.07f, -0.1f, -0.03f), pieL = V(-0.2f, 0, 0.06f), pieR = V(0.1f, 0, -0.08f), adelante = -10, lado = 16, giro = 8, cabeza = -16, cabezaGiro = -26, cejas = 0.8f, boca = 0.5f };
            p.L = Ir(-1, V(0.56f, 0.44f + late, 0.04f), V(0.4f, -1f, 0f), V(0.75f, 0.75f, 0.05f), V(-0.3f, 0.4f, -1f), Senala);
            p.R = Ir(1, V(-0.03f, 0.13f + late, 0.3f), V(1f, -0.25f, 0.1f), V(-0.8f, 0.72f, 0.05f), V(0.5f, 0.75f, -0.3f), Senala);
            return p;
        }

        // «Después se sienta»: en el pasto, con las piernas estiradas y apoyado atrás en las manos. Dura 3 s, con el levantarse.
        public const float SientaDura = 3f;
        public static PosePeon Sienta(float t)
        {
            float a = S(t / 0.45f) * (1 - S((t - 2.55f) / 0.45f)), mueve = Mathf.Sin(t * 5f);
            var p = new PosePeon
            {
                pies = 1, cadera = V(0, -0.86f * a, -0.12f * a), pieL = V(-0.05f, 0.03f * a, 0.76f * a), pieR = V(0.05f, (0.03f + 0.1f * Mathf.Sin(a * Mathf.PI)) * a, 0.8f * a), puntaL = (62 + 7 * mueve) * a, puntaR = (62 - 7 * mueve) * a,
                adelante = -20 * a + 30 * Mathf.Sin(a * Mathf.PI), cabeza = 8 * a, cejas = 0.3f, ojos = 0.35f * a,
            };
            for (int l = -1; l <= 1; l += 2)
            {
                var b = Ir(l, V(0.3f, -0.5f, -0.2f), V(0.5f, 0f, -1f), V(0.7f, -0.25f, -0.7f), V(0.6f, 0f, 0.7f), Abierta);
                b.usa = a;
                if (l < 0) p.L = b; else p.R = b;
            }
            return p;
        }

        // En el aire, saltando la valla.
        public static PosePeon Brinco()
        {
            var p = new PosePeon { adelante = 12, cabeza = -4 };
            for (int l = -1; l <= 1; l += 2)
            {
                var a = Ir(l, V(0.5f, -0.02f, 0.18f), V(0.4f, -1f, -0.4f), V(0.9f, 0.2f, 0.3f), V(0f, 0.6f, 1f), Abierta);
                a.usa = 0.8f;
                if (l < 0) p.L = a; else p.R = a;
            }
            return p;
        }
    }
}

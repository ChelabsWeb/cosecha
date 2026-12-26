// El caño de vacío (PROGRESION.md, tanda 4). Funciones puras: las usan el juego, la vista, el HUD y los tests.
// Se compra en el mostrador ($30.000, PROVISORIO) cuando abrís el cuarto corral (Cof Cof Frutilla). Desde ahí cada corral abierto tiene
// una boca con embudo contra la tranquera: le tirás con el clic derecho como a una tolva y el caño se lo lleva al club.
// El caño sube por un poste, cruza al medio del camino colgado de unos arcos a 3,4 m y baja a la tolva del club.
// Solo lo usás vos (y el dron): los empleados siguen descargando en las tolvas.
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha
{
    public static class Cano
    {
        public const string Item = "cano";
        public const float Costo = 30000;
        public const int DesdeCorral = 3;          // se vende cuando abrís Cof Cof Frutilla
        public const float Alto = 3.4f;            // a qué altura cruza el caño el camino
        public const float Radio = 0.075f;
        public const float Codo = 0.45f;           // radio de las curvas
        public const float Antes = 2.4f;           // a cuántos metros de la tolva del club dobla hacia ella
        public const float Caida = 1.0f;           // la punta queda a esto sobre la boca de la tolva
        public const float Velocidad = 28f;        // (15 hasta el 26/12: el caño pasó de 45 a 200 m) m/s del bulto que viaja por adentro
        public const float Pegados = 0.12f;        // tiros que entran más juntos que esto viajan en el mismo bulto

        public static bool Tiene(GameState s) => s != null && s.Has(Item);
        public static bool Vende(GameState s) => s != null && s.Plantas(DesdeCorral) > 0;
        // El corral c tiene boca andando: tenés el caño y el corral está abierto.
        public static bool Abierta(GameState s, int c) => Tiene(s) && s.Plantas(c) > 0;

        // Dónde va la boca: afuera de la valla, al costado del pórtico que no tiene el pizarrón (el cartel queda del lado del club).
        public static Vector2 Lugar(int c) => Corrales.Tranquera(c) + new Vector2(0.38f * Corrales.HaciaCamino(c), Corrales.Pilar + 0.9f);
        // La boca mira al club; el caño sube por detrás (del lado del fondo), sin meterse en el corral.
        public static Vector2 Frente(int c) => new Vector2(0, -1);

        // La boca andando más cercana, o -1.
        public static int Cercana(GameState s, Vector3 desde, IReadOnlyList<Vector3> bocas)
        {
            int best = -1; float bd = float.MaxValue;
            for (int c = 0; c < bocas.Count; c++)
            {
                if (!Abierta(s, c)) continue;
                float d = Plano(desde - bocas[c]);
                if (d < bd) { bd = d; best = c; }
            }
            return best;
        }

        // El corral abierto más lejano: hasta ahí llega el caño del medio del camino.
        public static int Ultimo(GameState s)
        {
            int u = -1;
            for (int c = 0; c < Razas.Count; c++) if (s != null && s.Plantas(c) > 0) u = c;
            return u;
        }

        // Dónde dobla hacia la tolva del club: un poco antes, para no pasar por arriba del mostrador.
        public static float ZCodo(Vector3 tolva) => tolva.z + Antes;

        // El caño del medio: de la punta (sobre la boca más lejana) al club, dobla hacia la tolva y baja.
        public static List<Vector3> Tronco(float zPunta, Vector3 tolva)
        {
            float zc = ZCodo(tolva);
            return new List<Vector3>
            {
                new Vector3(0, Alto, Mathf.Max(zPunta, zc + 1f)), new Vector3(0, Alto, zc), new Vector3(tolva.x, Alto, zc),
                new Vector3(tolva.x, Alto, tolva.z), new Vector3(tolva.x, tolva.y + Caida, tolva.z),
            };
        }

        // El ramal de una boca: sube de la salida del poste a la altura del caño y cruza hasta el medio del camino.
        public static List<Vector3> Ramal(Vector3 salida) => new List<Vector3>
        {
            salida, new Vector3(salida.x, Alto, salida.z), new Vector3(0, Alto, salida.z),
        };

        // Lo que recorre un tiro: el ramal y después el tronco desde donde entra el ramal hasta la tolva.
        public static List<Vector3> Ruta(Vector3 salida, Vector3 tolva)
        {
            var r = Ramal(salida);
            var t = Tronco(salida.z, tolva);
            for (int i = 1; i < t.Count; i++) r.Add(t[i]);
            return r;
        }

        // Los arcos que cuelgan el tronco: en los pasillos entre corrales que el caño cruza (x, z, giro en grados: 0 = los
        // postes a los lados del camino). El tramo que va a la tolva no lleva: un poste ahí tapa el mostrador.
        static readonly float[] Pasillos = ArmarPasillos();
        static float[] ArmarPasillos()
        {
            // uno antes del primer corral y cuatro en cada campo libre entre parcelas: el tramo más largo sin arco es el que
            // pasa por delante de un corral
            var z = new List<float> { Corrales.Arranque - 1.45f };
            float borde = (Corrales.Cada - Corrales.Largo) / 2 - 1.2f;
            for (int p = 0; p < Corrales.Huecos; p++)
                foreach (float d in new[] { -borde, -borde / 3, borde / 3, borde }) z.Add(Corrales.ZHueco(p) + d);
            return z.ToArray();
        }
        public const float AnchoArco = 1.65f;      // a cuánto del eje quedan los postes del modelo (Arco del caño)
        // El camino se ensanchó (25/12): el arco se estira a lo ancho para que los postes queden pasando las vallas.
        public static float EstiraArco => (Corrales.MedioCamino + 0.15f) / AnchoArco;
        public static List<Vector3> Arcos(float zPunta, Vector3 tolva)
        {
            var a = new List<Vector3>();
            float zc = ZCodo(tolva);
            foreach (var z in Pasillos) if (z > zc + 1f && z < zPunta - 0.5f) a.Add(new Vector3(0, z, 0));
            return a;
        }

        static float Plano(Vector3 d) => Mathf.Sqrt(d.x * d.x + d.z * d.z);
    }

    // Tubos por una polilínea: curvas redondeadas, el largo y el punto a cierta distancia del principio.
    public static class Tubo
    {
        // Cambia cada esquina por un arco de radio r (o lo que entre, si los tramos son cortos).
        public static List<Vector3> Redondear(IReadOnlyList<Vector3> p, float r, int pasos = 6)
        {
            var o = new List<Vector3>();
            if (p.Count == 0) return o;
            o.Add(p[0]);
            for (int i = 1; i < p.Count - 1; i++)
            {
                Vector3 a = p[i - 1], b = p[i], c = p[i + 1];
                Vector3 d0 = b - a, d1 = c - b;
                float l0 = d0.magnitude, l1 = d1.magnitude;
                if (l0 < 1e-4f || l1 < 1e-4f) continue;
                d0 /= l0; d1 /= l1;
                float cos = Mathf.Clamp(Vector3.Dot(d0, d1), -1f, 1f);
                if (cos > 0.9995f) { o.Add(b); continue; }
                float k = Mathf.Min(r, l0 * 0.49f, l1 * 0.49f);
                Vector3 e0 = b - d0 * k, e1 = b + d1 * k;
                for (int s = 0; s <= pasos; s++)
                {
                    float t = s / (float)pasos;
                    // Bézier cuadrática con la esquina de control: sale tangente a los dos tramos
                    o.Add((1 - t) * (1 - t) * e0 + 2 * (1 - t) * t * b + t * t * e1);
                }
            }
            if (p.Count > 1) o.Add(p[p.Count - 1]);
            return o;
        }

        public static float Largo(IReadOnlyList<Vector3> p)
        {
            float l = 0;
            for (int i = 1; i < p.Count; i++) l += Vector3.Distance(p[i - 1], p[i]);
            return l;
        }

        // El punto a s metros del principio (y hacia dónde va el tubo ahí).
        public static Vector3 En(IReadOnlyList<Vector3> p, float s, out Vector3 dir)
        {
            dir = Vector3.forward;
            if (p.Count == 0) return Vector3.zero;
            if (p.Count == 1 || s <= 0) { if (p.Count > 1) dir = (p[1] - p[0]).normalized; return p[0]; }
            for (int i = 1; i < p.Count; i++)
            {
                float l = Vector3.Distance(p[i - 1], p[i]);
                if (l < 1e-6f) continue;
                dir = (p[i] - p[i - 1]) / l;
                if (s <= l) return p[i - 1] + dir * s;
                s -= l;
            }
            return p[p.Count - 1];
        }

        // Malla de un tubo por la polilínea (ya redondeada). Marcos que viajan sin torcerse; tapas planas si se piden.
        public static void Malla(IReadOnlyList<Vector3> p, float r, int lados, List<Vector3> v, List<Vector3> n, List<int> tri,
                                 bool tapa0 = false, bool tapa1 = false)
        {
            if (p.Count < 2) return;
            Vector3 t0 = (p[1] - p[0]).normalized;
            Vector3 u = Vector3.Cross(t0, Mathf.Abs(t0.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            int base0 = v.Count;
            for (int i = 0; i < p.Count; i++)
            {
                Vector3 ta = i > 0 ? (p[i] - p[i - 1]).normalized : t0;
                Vector3 tb = i < p.Count - 1 ? (p[i + 1] - p[i]).normalized : ta;
                Vector3 t = (ta + tb).normalized; if (t.sqrMagnitude < 1e-6f) t = tb;
                u = (u - Vector3.Dot(u, t) * t).normalized;
                Vector3 w = Vector3.Cross(t, u);
                // en una curva el anillo se estira para que el caño no se afine
                float k = 1f / Mathf.Max(0.5f, Vector3.Dot(ta, t));
                for (int j = 0; j <= lados; j++)
                {
                    float a = j / (float)lados * Mathf.PI * 2;
                    Vector3 d = u * Mathf.Cos(a) + w * Mathf.Sin(a);
                    v.Add(p[i] + d * (r * Escala(d, ta, tb, k)));
                    n.Add(d);
                }
            }
            int fila = lados + 1;
            for (int i = 0; i < p.Count - 1; i++)
                for (int j = 0; j < lados; j++)
                {
                    int a = base0 + i * fila + j, b = a + fila;
                    tri.Add(a); tri.Add(b); tri.Add(a + 1);
                    tri.Add(a + 1); tri.Add(b); tri.Add(b + 1);
                }
            if (tapa0) Tapa(p[0], -(p[1] - p[0]).normalized, base0, fila, lados, v, n, tri, true);
            if (tapa1) Tapa(p[p.Count - 1], (p[p.Count - 1] - p[p.Count - 2]).normalized, base0 + (p.Count - 1) * fila, fila, lados, v, n, tri, false);
        }

        // En las curvas el anillo va inclinado (sigue la bisectriz): se estira en el plano de la curva para no estrangular el caño.
        static float Escala(Vector3 d, Vector3 ta, Vector3 tb, float k)
        {
            Vector3 eje = tb - ta;
            if (eje.sqrMagnitude < 1e-6f) return 1f;
            eje.Normalize();
            float c = Mathf.Abs(Vector3.Dot(d, eje));
            return Mathf.Lerp(1f, k, c);
        }

        static void Tapa(Vector3 c, Vector3 afuera, int anillo, int fila, int lados, List<Vector3> v, List<Vector3> n, List<int> tri, bool inicio)
        {
            int ci = v.Count;
            v.Add(c); n.Add(afuera);
            int b = v.Count;
            for (int j = 0; j <= lados; j++) { v.Add(v[anillo + j]); n.Add(afuera); }
            for (int j = 0; j < lados; j++)
            {
                if (inicio) { tri.Add(ci); tri.Add(b + j); tri.Add(b + j + 1); }
                else { tri.Add(ci); tri.Add(b + j + 1); tri.Add(b + j); }
            }
        }
    }
}

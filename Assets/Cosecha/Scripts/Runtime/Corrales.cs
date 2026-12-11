// Dónde va cada corral: dos columnas a los lados del camino que sale del club, de a pares, cada par más lejos de la tolva.
// Coordenadas en planta (x, z) de Unity. Función pura: la usan el editor (terreno, vallas) y el juego (plantas, cartel).
using UnityEngine;

namespace Cosecha
{
    public static class Corrales
    {
        public static readonly Vector2 Tolva = new Vector2(0, -8.45f);
        public const float Paso = 1.4f, Margen = 0.9f;                 // entre plantas · de la última planta a la valla
        public const int PorFila = 4;
        public const float Lado = (PorFila - 1) * Paso + 2 * Margen;    // 6 m
        static readonly Vector2[] Centro =
        {
            new Vector2(-4.5f, 3.2f), new Vector2(4.5f, 3.2f),
            new Vector2(-4.5f, 11.1f), new Vector2(4.5f, 11.1f),
            new Vector2(-4.5f, 19.0f), new Vector2(4.5f, 19.0f),
        };

        public static Vector2 CentroDe(int c) => Centro[c];
        public static Rect Valla(int c) => new Rect(Centro[c] - Vector2.one * (Lado / 2), Vector2.one * Lado);
        public static float DistanciaTolva(int c) => Vector2.Distance(Centro[c], Tolva);

        // La planta k (0..15): fila por fila, empezando por la más cercana a la tolva.
        public static Vector2 Planta(int c, int k)
        {
            int fila = k / PorFila, col = k % PorFila;
            return Centro[c] + new Vector2((col - (PorFila - 1) * 0.5f) * Paso, (fila - (PorFila - 1) * 0.5f) * Paso);
        }

        // 1 hacia el camino central, -1 hacia afuera
        public static float HaciaCamino(int c) => Centro[c].x < 0 ? 1 : -1;

        // Centro de la tranquera, sobre la valla que da al camino.
        public static Vector2 Tranquera(int c)
        {
            var r = Valla(c);
            return new Vector2(Centro[c].x < 0 ? r.xMax : r.xMin, Centro[c].y);
        }

        // El cartel: afuera, al costado de la tranquera, del lado de la tolva.
        public static Vector2 Cartel(int c) => Tranquera(c) + new Vector2(0.55f * HaciaCamino(c), -1.7f);

        // Hacia dónde mira la cara del cartel: al camino. Así la tabla queda paralela a la valla.
        public static Vector2 CartelFrente(int c) => new Vector2(HaciaCamino(c), 0);

        // El cartel al alcance que el jugador está mirando (los de cada par quedan enfrentados a 1,9 m),
        // o -1. Manda la dirección; la distancia solo desempata.
        public static int CartelMirado(Vector2 pos, Vector2 mira, float alcance)
        {
            int best = -1; float bs = float.NegativeInfinity;
            for (int c = 0; c < Centro.Length; c++)
            {
                var d = Cartel(c) - pos; float m = d.magnitude;
                if (m >= alcance) continue;
                float s = (m > 1e-4f ? Vector2.Dot(mira, d / m) : 1f) - 0.15f * m;
                if (s > bs) { bs = s; best = c; }
            }
            return best;
        }

        // Índice del corral que contiene el punto, o -1.
        public static int En(Vector2 p, float pad = 0)
        {
            for (int c = 0; c < Centro.Length; c++)
            {
                var r = Valla(c);
                if (p.x > r.xMin - pad && p.x < r.xMax + pad && p.y > r.yMin - pad && p.y < r.yMax + pad) return c;
            }
            return -1;
        }

        // Rectángulo que abarca todos los corrales.
        public static Rect Todo
        {
            get
            {
                var r = Valla(0);
                for (int c = 1; c < Centro.Length; c++) { var v = Valla(c); r = Rect.MinMaxRect(Mathf.Min(r.xMin, v.xMin), Mathf.Min(r.yMin, v.yMin), Mathf.Max(r.xMax, v.xMax), Mathf.Max(r.yMax, v.yMax)); }
                return r;
            }
        }
    }
}

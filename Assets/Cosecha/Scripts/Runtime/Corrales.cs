// Dónde va cada corral: uno a cada lado del camino que sale del club, de a uno, cada parcela más lejos que la anterior.
// 26/12 (ROADMAP §9): antes iban de a pares y pegados; ahora hay 36 m de una parcela a la otra. El primero no se movió.
// Coordenadas en planta (x, z) de Unity. Función pura: la usan el editor (terreno, vallas) y el juego (plantas, cartel).
using UnityEngine;

namespace Cosecha
{
    public static class Corrales
    {
        public static readonly Vector2 Tolva = new Vector2(0, -8.45f);
        // 25/12, pedido del usuario: «corrales mucho más grandes, muchísimas más plantas». Cada corral pasa de 4×4 (16 plantas,
        // 6 m de lado) a PorFila × Filas. 26/12, con el mapa grande: «los corrales tienen que ser más grandes entonces»: de 8 × 8
        // (10,9 m) a 16 × 16 (21,3 m), cuatro veces la superficie. Se compran de a dos surcos enteros (Economy.Compra).
        public const float Paso = 1.3f, Margen = 0.9f;                 // entre plantas · de la última planta a la valla
        public const int PorFila = 16;                                  // plantas por surco (a lo ancho, en x)
        public const int Filas = 16;                                    // surcos por corral (a lo largo, en z)
        public const int Plantas = PorFila * Filas;                     // 256
        public const float Ancho = (PorFila - 1) * Paso + 2 * Margen;   // 21,3 m en x
        public const float Largo = (Filas - 1) * Paso + 2 * Margen;     // 21,3 m en z
        public const float MedioCamino = 2.0f;                          // del eje del camino a la valla de cada lado
        public const float Cada = 36f;                                  // de una parcela a la siguiente, a lo largo del camino
        public const float Arranque = 0.4f;                             // z de la primera valla, la que mira al club
        public const float Hueco = 3.2f;                                // ancho libre de la entrada (el portón de dos hojas)
        public const float Pilar = Hueco / 2 + 0.25f;                   // del medio de la entrada al eje de cada pilar del pórtico
        public const int Cuantos = 6, Huecos = Cuantos - 1;
        public const float ZFondo = Arranque + Huecos * Cada + Largo;   // z de la última valla (201,7)
        static readonly Vector2[] Centro = Centros();

        static Vector2[] Centros()
        {
            var c = new Vector2[Cuantos];
            for (int i = 0; i < c.Length; i++)
                c[i] = new Vector2((i % 2 == 0 ? -1 : 1) * (MedioCamino + Ancho / 2), Arranque + Largo / 2 + i * Cada);
            return c;
        }

        public static Vector2 CentroDe(int c) => Centro[c];
        public static Rect Valla(int c) => new Rect(Centro[c] - new Vector2(Ancho, Largo) / 2, new Vector2(Ancho, Largo));
        public static float DistanciaTolva(int c) => Vector2.Distance(Centro[c], Tolva);
        // El medio del campo libre que queda entre la parcela p y la siguiente.
        public static float ZHueco(int p) => Arranque + Largo / 2 + (p + 0.5f) * Cada;

        // La planta k (0..Plantas-1): surco por surco, empezando por el más cercano a la tolva.
        public static Vector2 Planta(int c, int k)
        {
            int fila = k / PorFila, col = k % PorFila;
            return Centro[c] + new Vector2((col - (PorFila - 1) * 0.5f) * Paso, (fila - (Filas - 1) * 0.5f) * Paso);
        }

        // 1 hacia el camino central, -1 hacia afuera
        public static float HaciaCamino(int c) => Centro[c].x < 0 ? 1 : -1;

        // Centro de la tranquera, sobre la valla que da al camino.
        public static Vector2 Tranquera(int c)
        {
            var r = Valla(c);
            return new Vector2(Centro[c].x < 0 ? r.xMax : r.xMin, Centro[c].y);
        }

        // El pizarrón: afuera, al costado del pórtico, del lado de la tolva.
        public static Vector2 Cartel(int c) => Tranquera(c) + new Vector2(0.55f * HaciaCamino(c), -(Pilar + 1.2f));

        // Hacia dónde mira la cara del cartel: al camino. Así la tabla queda paralela a la valla.
        public static Vector2 CartelFrente(int c) => new Vector2(HaciaCamino(c), 0);

        // El cartel al alcance que el jugador está mirando, o -1. Manda la dirección; la distancia solo desempata.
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

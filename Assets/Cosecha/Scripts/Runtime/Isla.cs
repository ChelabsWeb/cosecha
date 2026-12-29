// La isla (ROADMAP §9.6, punto 3, 28/12): todo lo que hay del alambrado para afuera. La franja de juego no cambia.
// Al este y al sur, playa y mar abierto; al oeste, una loma verde; al norte, el volcán (Paisaje.AlturaCerro). Al suroeste,
// la caleta: una playa a la que se puede ir, con el muelle, el sendero desde el club y el lote para la casa.
// Dónde está la costa, qué altura tiene, hasta dónde se camina y qué islas se ven a lo lejos. Funciones puras: las usan el
// terreno (GroundShape), el armado de la escena (SceneBuilder.Isla.cs), el juego y los tests.
using UnityEngine;

namespace Cosecha
{
    public static class Isla
    {
        // ---------- la costa ----------
        public const float Mar = -1.5f;                 // el nivel del agua (el suelo de la chacra está en 0)
        public const float Playa = 13f;                 // metros de arena, de la orilla al pasto
        public const float CostaMar = 52f;              // del eje del camino a la orilla, del lado del mar abierto
        public const float CostaLoma = 106f;            // y del lado de la loma
        public const float CostaVaria = 5f, CostaPuntas = 15f;   // cuánto entra (bahías) y cuánto sale (puntas) la orilla
        public const float HondoMax = 5f;               // hasta dónde baja el fondo

        // Cuánto manda la loma en ese lado (0 = mar abierto, 1 = loma): al oeste, del tajamar para el norte.
        public static float Loma(float x, float z) => Paisaje.Escalon(10f, -22f, x) * Paisaje.Escalon(0f, 44f, z);

        // Metros tierra adentro desde la orilla (negativo: en el agua). Adentro del alambrado siempre da más que la playa.
        public static float Tierra(float x, float z)
        {
            float calma = Paisaje.Escalon(16f, 36f, Vector2.Distance(new Vector2(x, z), Caleta));   // en la caleta la orilla es pareja
            float n = (GroundShape.Fbm(x * 0.035f + 60, z * 0.035f - 20, 3) - 0.4375f) * 2.6f;
            float d = Mathf.Lerp(CostaMar, CostaLoma, Loma(x, z)) + n * (n > 0 ? CostaPuntas : CostaVaria) * calma - GroundShape.Radio(x, z);
            // el volcán trae su propia costa: la que sea mayor, empalmadas con una curva
            float v = Paisaje.CerroAncho + 15f + n * 3f - Vector2.Distance(new Vector2(x, z), Paisaje.Cerro);
            const float k = 14f; float h = Mathf.Max(k - Mathf.Abs(d - v), 0) / k;
            return Mathf.Max(d, v) + h * h * k * 0.25f;
        }

        // La altura del terreno cerca del agua: recibe la de tierra firme y la empalma con la playa y el fondo del mar.
        public static float Altura(float h, float d)
        {
            if (d >= Playa) return h;
            if (d <= 0) return Mar - HondoMax * (1 - Mathf.Exp(d * 0.13f / HondoMax * 1.6f));
            float t = d / Playa, arena = Mar * (1 - t) * (1 - t * 0.35f);
            return Mathf.Lerp(arena, h, Paisaje.Escalon(0.4f, 1f, t));
        }

        // Cuánta arena hay (0..1), con el borde del pasto comido.
        public static float Arena(float x, float z)
        {
            if (GroundShape.Radio(x, z) < GroundShape.PlayR - 6f) return 0;
            float n = GroundShape.Fbm(x * 0.35f + 12, z * 0.35f - 6, 3) - 0.44f;
            return 1 - Paisaje.Escalon(Playa * 0.62f, Playa * 0.92f, Tierra(x, z) + n * 7f);
        }

        // ---------- la caleta ----------
        // El sendero sale de la explanada del club, pasa el alambrado y termina en el muelle.
        public static readonly Vector2[] Sendero = { new Vector2(-6.6f, -6.6f), new Vector2(-18f, -4.6f), new Vector2(-29f, -6.8f), new Vector2(-41.5f, -6f) };
        public const float SenderoMedio = 0.95f;
        public static readonly Vector2 MuelleDesde = new Vector2(-41f, -6f), MuelleHasta = new Vector2(-61f, -6f);
        public const float MuelleMedio = 1.15f, MuelleAlto = -0.55f;    // la mitad del ancho y la altura de las tablas
        public static readonly Vector2 Caleta = new Vector2(-46f, -7f);
        public static readonly Vector2 Lote = new Vector2(-31.5f, -14.5f);  // donde va la casa (punto 5 de las ideas del 28/12)
        public const float LoteR = 6f;

        public static float AlSendero(Vector2 p)
        {
            float m = float.MaxValue;
            for (int i = 0; i + 1 < Sendero.Length; i++) m = Mathf.Min(m, AlTramo(p, Sendero[i], Sendero[i + 1], out _));
            return m;
        }
        static float AlTramo(Vector2 p, Vector2 a, Vector2 b, out Vector2 q)
        {
            Vector2 d = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude);
            q = a + d * t; return Vector2.Distance(p, q);
        }

        // ---------- hasta dónde se camina ----------
        // La franja de juego y, pegadas, las partes de la caleta: el paso del alambrado, la orilla, el lote y el muelle. Cada
        // una es un tramo con un radio; estás afuera si no estás en ninguna.
        struct Parte { public Vector2 a, b; public float r; public bool muelle; }
        static readonly Parte[] Partes =
        {
            new Parte { a = GroundShape.PlayC, b = GroundShape.Norte, r = GroundShape.PlayLim },
            new Parte { a = new Vector2(-24f, -6f), b = new Vector2(-29f, -6.8f), r = 1.9f },
            new Parte { a = new Vector2(-29f, -6.8f), b = new Vector2(-42f, -6f), r = 1.9f },
            new Parte { a = new Vector2(-39.5f, -16f), b = new Vector2(-45f, 3f), r = 5.2f },
            new Parte { a = Lote, b = new Vector2(-39f, -9f), r = LoteR },
            new Parte { a = MuelleDesde, b = MuelleHasta, r = MuelleMedio - 0.3f, muelle = true },
        };

        // Cuántos metros afuera de lo caminable está (negativo: adentro) y el lugar permitido más cercano. margen achica todo.
        public static float Afuera(Vector2 p, out Vector2 adentro, float margen = 0, bool rodando = false)
        {
            float mejor = float.MaxValue; adentro = p;
            foreach (var k in Partes)
            {
                if (k.muelle && rodando) continue;                 // con ruedas, al muelle no
                float d = AlTramo(p, k.a, k.b, out var q) - Mathf.Max(0.05f, k.r - margen);
                if (d >= mejor) continue;
                mejor = d; adentro = d <= 0 ? p : p + (q - p).normalized * d;
                if (d <= 0) return d;
            }
            return mejor;
        }
        public static bool Adentro(Vector2 p, float margen = 0) => Afuera(p, out _, margen) <= 0;
        // ¿Está en la caleta (del otro lado del alambrado)?
        public static bool EnCaleta(Vector2 p) => GroundShape.Radio(p.x, p.y) > GroundShape.PlayLim + 0.05f && p.x < 0 && p.y < 12f && Adentro(p, -0.3f);
        // ¿Está arriba de las tablas del muelle?
        public static bool EnMuelle(Vector2 p) => p.x < MuelleDesde.x && p.x > MuelleHasta.x - MuelleMedio && Mathf.Abs(p.y - MuelleDesde.y) <= MuelleMedio;
        // ¿El alambrado se corta acá para dejar pasar el sendero?
        public const float PasoMedio = 1.7f;
        public static bool EnElPaso(Vector2 p) => p.x < 0 && AlTramo(p, Sendero[1], Sendero[2], out _) < PasoMedio;
        // ¿Hay que dejarlo libre de monte? El sendero, el lote, la playa que se camina y la vista del muelle.
        public static bool Despejado(Vector2 p, float pad) => p.x < -6 && p.y < 14 && (AlSendero(p) < SenderoMedio + pad || Vector2.Distance(p, Lote) < LoteR + pad || AlTramo(p, Partes[3].a, Partes[3].b, out _) < Partes[3].r + pad);

        // ---------- las islas del horizonte ----------
        public struct Vecina { public Vector2 en; public float ancho, alto, giro; }
        public static readonly Vecina[] Vecinas =
        {
            new Vecina { en = new Vector2(262f, 150f), ancho = 58f, alto = 30f, giro = 20f },
            new Vecina { en = new Vector2(318f, 96f), ancho = 34f, alto = 15f, giro = -15f },
            new Vecina { en = new Vector2(205f, -165f), ancho = 72f, alto = 38f, giro = 50f },
            new Vecina { en = new Vector2(-70f, -330f), ancho = 46f, alto = 20f, giro = 5f },
            new Vecina { en = new Vector2(30f, -372f), ancho = 80f, alto = 44f, giro = -8f },
            new Vecina { en = new Vector2(-318f, -120f), ancho = 60f, alto = 27f, giro = 80f },
        };
        // El perfil de una isla lejana: k va de 0 (el centro) a 1 (la orilla) y a es el rumbo. De 0 a 1.
        public static float PerfilVecina(int i, float k, float a)
        {
            float n = GroundShape.Noise(Mathf.Cos(a) * 2.1f + i * 7.7f, Mathf.Sin(a) * 2.1f + i * 3.1f);
            float loma = Mathf.Pow(Mathf.Clamp01(1 - k), 1.25f) * (0.72f + 0.5f * n);
            float punta = 0.55f * Mathf.Exp(-Mathf.Pow((k - 0.45f) / 0.16f, 2)) * Paisaje.Escalon(0.55f, 0.8f, n);   // un segundo cerro, al costado
            return Mathf.Clamp01(loma + punta);
        }
    }
}
